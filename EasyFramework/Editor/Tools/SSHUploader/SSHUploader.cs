using UnityEditor;

namespace EasyFramework.Editor
{
    public class SSHUploader : ToolBase<SSHUploader>
    {
        private bool _synchronous;

        public override int Order => ToolOrder.SSHUploader;

        protected override void OnSelfExecute()
        {
            if (_synchronous) SSHUploaderUtility.UploadSync(SSHUploaderSettings.Instance);
            else SSHUploaderUtility.Upload(SSHUploaderSettings.Instance);
        }

        public void ExecuteSync()
        {
            _synchronous = true;
            try { Execute(); }
            finally { _synchronous = false; }
        }

        [MenuItem("EasyFramework/Tools/SSHUploader - Execute", priority = ToolOrder.SSHUploader)]
        public static void MenuItem() => Instance.Execute();

        [MenuItem("EasyFramework/Tools/SSHUploader - Execute Sync", priority = ToolOrder.SSHUploader + 1)]
        public static void MenuItemSync() => Instance.ExecuteSync();
    }
}
