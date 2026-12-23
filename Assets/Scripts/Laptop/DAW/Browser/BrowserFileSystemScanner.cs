using UnityEngine;
using System.IO;
using System;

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
        string[] subDirectories;
        string[] files;
        try
        {
            subDirectories = Directory.GetDirectories(parentNode.FullPath);
            files = Directory.GetFiles(parentNode.FullPath);
        }
        catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
        {
            Debug.LogWarning($"Cannot read sample folder {parentNode.FullPath}: {exception.Message}");
            return;
        }
        foreach (string dirPath in subDirectories)
        { 
            try
            {
                if ((File.GetAttributes(dirPath) & FileAttributes.ReparsePoint) != 0) continue;
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                continue;
            }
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
