using System.Collections.Generic;
using UnityEngine;

// Class này đại diện cho một từ khóa trên bảng
[System.Serializable]
public class WordData
{
    public string word;       // Từ khóa (VD: "ANI")
    public int startX;        // Tọa độ X trên lưới
    public int startY;        // Tọa độ Y trên lưới
    public bool isVertical;   // True nếu đặt dọc, False nếu đặt ngang
}

// Class này đại diện cho toàn bộ dữ liệu của một màn chơi
[System.Serializable]
public class LevelData
{
    public string levelLetters;       // Các chữ cái ở vòng tròn dưới (VD: "A,I,N")
    public List<WordData> words;      // Danh sách các từ cần ghép
}

// --- THÊM CLASS NÀY ĐỂ UNITY ĐỌC ĐƯỢC FILE JSON ---
[System.Serializable]
public class LevelCollection
{
    public List<LevelData> levels;
}