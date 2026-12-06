using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class WordData
{
    public string word;
    public string meaning;
    public int startX;
    public int startY;
    public bool isVertical;
}

[System.Serializable]
public class LevelData
{
    public string levelLetters;
    public string topic;
    public string mode;
    public int timeLimit;
    public List<WordData> words;
}

[System.Serializable]
public class LevelCollection
{
    public List<LevelData> levels;
}