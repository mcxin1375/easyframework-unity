using System;

namespace EasyFramework.Tests
{
    [ProjectSettings(ProjectSettingsAttribute.ETag.Editor)]
    public sealed class ProjectSettingsEditorFixture : ProjectSettings<ProjectSettingsEditorFixture>
    {
        public int value = 7;
        [NonSerialized] public int onCreateCount;

        protected override void OnCreate() => onCreateCount++;
    }
}
