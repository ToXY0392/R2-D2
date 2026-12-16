using Microsoft.VisualBasic.FileIO;

namespace R2.Core;

public interface IRecycleBin
{
    void Send(string path);
}

public sealed class WindowsRecycleBin : IRecycleBin
{
    public void Send(string path)
    {
        // USB sticks and network drives have no Recycle Bin: deleting there would be final, so it is refused.
        if (new DriveInfo(Path.GetPathRoot(path)!).DriveType != DriveType.Fixed)
            throw new FileRefusedException("Ce lecteur n’a pas de Corbeille : la suppression serait définitive.");
        if (Directory.Exists(path)) FileSystem.DeleteDirectory(path, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
        else FileSystem.DeleteFile(path, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
    }
}
