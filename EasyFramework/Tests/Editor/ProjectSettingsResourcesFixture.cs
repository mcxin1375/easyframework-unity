using System;

namespace EasyFramework.Tests
{
    [ProjectSettings(ProjectSettingsAttribute.ETag.Resources)]
    public sealed class ProjectSettingsResourcesFixture : ProjectSettings<ProjectSettingsResourcesFixture>
    {
        public int value;
        [NonSerialized] public int onCreateCount;

        protected override void OnCreate() => onCreateCount++;
    }
}
