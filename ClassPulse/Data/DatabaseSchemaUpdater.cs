using At.luki0606.ClassPulse.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.EntityFrameworkCore.Storage;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Globalization;

namespace At.luki0606.ClassPulse.Data
{
    /// <summary>
    /// Brings an existing SQLite database in line with the current EF model.
    /// <see cref="Microsoft.EntityFrameworkCore.Infrastructure.DatabaseFacade.EnsureCreated"/> only creates a database that does not exist yet,
    /// so columns added to entities later would be missing in existing databases.
    /// This adds every missing column (additive changes only - no renames or removals).
    /// </summary>
    public static class DatabaseSchemaUpdater
    {
        private static readonly Guid _mathSubjectId = Guid.Parse("00000000-0000-0000-0000-000000000001");
        private static readonly Guid _germanSubjectId = Guid.Parse("00000000-0000-0000-0000-000000000002");
        private static readonly Guid _generalStudiesSubjectId = Guid.Parse("00000000-0000-0000-0000-000000000003");

        /// <summary>
        /// Creates the database if it does not exist, seeds the default subjects for a newly created database in the active language,
        /// and then adds any missing columns.
        /// </summary>
        /// <param name="dbContext">The context of the database to update.</param>
        /// <param name="culture">The language used to seed default subjects for a newly created database, or <see langword="null"/> to use the active UI culture.</param>
        public static void EnsureCreatedAndUpToDate(AppDbContext dbContext, CultureInfo? culture = null)
        {
            if (dbContext.Database.EnsureCreated())
            {
                SeedDefaultSubjects(dbContext, culture);
            }

            AddMissingColumns(dbContext);
        }

        private static void SeedDefaultSubjects(AppDbContext dbContext, CultureInfo? culture)
        {
            CultureInfo effectiveCulture = culture ?? Resources.Resources.Culture ?? CultureInfo.CurrentUICulture;

            dbContext.Subjects.AddRange(
                new Subject(_mathSubjectId, GetSeedText("Seed_Subject_Math_Name", effectiveCulture), GetSeedText("Seed_Subject_Math_Code", effectiveCulture)),
                new Subject(_germanSubjectId, GetSeedText("Seed_Subject_German_Name", effectiveCulture), GetSeedText("Seed_Subject_German_Code", effectiveCulture)),
                new Subject(_generalStudiesSubjectId, GetSeedText("Seed_Subject_GeneralStudies_Name", effectiveCulture), GetSeedText("Seed_Subject_GeneralStudies_Code", effectiveCulture)));
            dbContext.SaveChanges();
        }

        private static string GetSeedText(string key, CultureInfo culture)
        {
            return Resources.Resources.ResourceManager.GetString(key, culture)
                ?? throw new InvalidOperationException($"Missing resource '{key}'.");
        }

        /// <summary>
        /// Adds every column of the EF model that is missing from an existing table. Missing tables are skipped.
        /// </summary>
        /// <param name="dbContext">The context of the database to update.</param>
        public static void AddMissingColumns(AppDbContext dbContext)
        {
            IMigrationsSqlGenerator sqlGenerator = dbContext.GetService<IMigrationsSqlGenerator>();
            IMigrationCommandExecutor commandExecutor = dbContext.GetService<IMigrationCommandExecutor>();
            IRelationalConnection relationalConnection = dbContext.GetService<IRelationalConnection>();

            DbConnection connection = dbContext.Database.GetDbConnection();
            bool openedHere = connection.State != ConnectionState.Open;
            if (openedHere)
            {
                connection.Open();
            }

            try
            {
                foreach (IEntityType entityType in dbContext.Model.GetEntityTypes())
                {
                    string? tableName = entityType.GetTableName();
                    if (tableName is null)
                    {
                        continue;
                    }

                    HashSet<string> existingColumns = GetExistingColumns(connection, tableName);
                    if (existingColumns.Count == 0)
                    {
                        // Table does not exist at all - not handled here.
                        continue;
                    }

                    StoreObjectIdentifier table = StoreObjectIdentifier.Table(tableName, entityType.GetSchema());

                    foreach (IProperty property in entityType.GetProperties())
                    {
                        string? columnName = property.GetColumnName(table);
                        if (columnName is null || existingColumns.Contains(columnName))
                        {
                            continue;
                        }

                        AddColumnOperation operation = BuildAddColumnOperation(entityType, tableName, property, columnName);
                        IReadOnlyList<MigrationCommand> commands = sqlGenerator.Generate([operation], dbContext.Model);
                        commandExecutor.ExecuteNonQuery(commands, relationalConnection);
                        existingColumns.Add(columnName);
                    }
                }
            }
            finally
            {
                if (openedHere)
                {
                    connection.Close();
                }
            }
        }

        private static HashSet<string> GetExistingColumns(DbConnection connection, string tableName)
        {
            HashSet<string> columns = new(StringComparer.OrdinalIgnoreCase);

            using DbCommand command = connection.CreateCommand();
            command.CommandText = "SELECT name FROM pragma_table_info(@tableName);";
            DbParameter parameter = command.CreateParameter();
            parameter.ParameterName = "@tableName";
            parameter.Value = tableName;
            command.Parameters.Add(parameter);

            using DbDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                columns.Add(reader.GetString(reader.GetOrdinal("name")));
            }

            return columns;
        }

        private static AddColumnOperation BuildAddColumnOperation(
            IEntityType entityType,
            string tableName,
            IProperty property,
            string columnName)
        {
            RelationalTypeMapping typeMapping = property.GetRelationalTypeMapping();
            string? defaultSql = property.GetDefaultValueSql();
            object? defaultValue = property.GetDefaultValue();

            if (defaultSql is null && defaultValue is null && !property.IsNullable)
            {
                // SQLite requires a default for NOT NULL columns added to existing tables.
                defaultValue = GetClrDefault(property.ClrType);
            }

            return new AddColumnOperation
            {
                Table = tableName,
                Schema = entityType.GetSchema(),
                Name = columnName,
                ClrType = Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType,
                ColumnType = property.GetColumnType() ?? typeMapping.StoreType,
                IsNullable = property.IsNullable,
                DefaultValueSql = defaultSql,
                DefaultValue = defaultValue
            };
        }

        private static object GetClrDefault(Type clrType)
        {
            Type type = Nullable.GetUnderlyingType(clrType) ?? clrType;
            if (type == typeof(string))
            {
                return string.Empty;
            }

            return Activator.CreateInstance(type)
                ?? throw new InvalidOperationException($"Cannot determine default value for {clrType}.");
        }
    }
}
