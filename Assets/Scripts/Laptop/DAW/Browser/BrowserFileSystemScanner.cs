using UnityEngine;
using System.IO;

public static class BrowserFileSystemScanner
{
    public static BrowserNode ScanDirectory(string rootPath)
    {
        if (!Directory.Exists(rootPath)) 
        {
            Debug.LogError($"Папка не найдена: {rootPath}");
            return null;
        }

        BrowserNode rootNode = new BrowserNode("Library", rootPath, BrowserNodeType.Folder);
        PopulateNode(rootNode);

        return rootNode;
    }

    private static void PopulateNode(BrowserNode parentNode)
    {
        string[] subDirectories = Directory.GetDirectories(parentNode.FullPath);
        foreach (string dirPath in subDirectories)
        { 
            string dirName = Path.GetFileName(dirPath);

            if (dirName.Contains("???") || dirName.Contains("LOCKED"))
            {
                BrowserNode lockedFolder = new BrowserNode(dirName, dirPath, BrowserNodeType.LockedFolder);
                // Заблокированная папка по сюжету
                lockedFolder.IsLocked = true;
                // 
                lockedFolder.LockDescription = "I/O ERROR: USB-порт поврежден. Требуется ремонт";
                parentNode.Children.Add(lockedFolder);
                continue;
            }

            BrowserNode folderNode = new BrowserNode(dirName, dirPath, BrowserNodeType.Folder);

            parentNode.Children.Add(folderNode);

            PopulateNode(folderNode);
        }

        string[] files = Directory.GetFiles(parentNode.FullPath);
        foreach (string filepath in files)
        {
            string extention = Path.GetExtension(filepath).ToLower(); 
            if (extention == ".wav" || extention == ".mp3")
            {
                // имя без расширения 
                string fileName = Path.GetFileNameWithoutExtension(filepath);

                BrowserNode audioNode = new BrowserNode(fileName, filepath, BrowserNodeType.AudioFile);

                parentNode.Children.Add(audioNode);
            }
        }
    }
}
