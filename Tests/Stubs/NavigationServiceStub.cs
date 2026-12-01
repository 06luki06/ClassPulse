using At.luki0606.ClassPulse.Services;
using At.luki0606.ClassPulse.ViewModels;

namespace At.luki0606.ClassPulse.Tests.Stubs
{
    internal sealed class NavigationServiceStub : INavigationService
    {
        public int HomeNavigationCount { get; private set; }

        public int SettingsNavigationCount { get; private set; }

        public List<ClassDetailViewModel> ClassDetailNavigations { get; } = [];

        public List<StudentDetailViewModel> StudentDetailNavigations { get; } = [];

        public void NavigateToHome()
        {
            HomeNavigationCount++;
        }

        public void NavigateToSettings()
        {
            SettingsNavigationCount++;
        }

        public void NavigateToClassDetail(ClassDetailViewModel classDetailViewModel)
        {
            ClassDetailNavigations.Add(classDetailViewModel);
        }

        public void NavigateToStudentDetail(StudentDetailViewModel studentDetailViewModel)
        {
            StudentDetailNavigations.Add(studentDetailViewModel);
        }
    }
}
