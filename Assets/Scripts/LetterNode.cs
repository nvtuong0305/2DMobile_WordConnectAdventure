using UnityEngine;
using UnityEngine.EventSystems;

public class LetterNode : MonoBehaviour, IPointerDownHandler, IPointerEnterHandler, IPointerUpHandler
{
    public char myLetter;
    private InputController controller;

    public void Setup(char letter, InputController ctrl)
    {
        myLetter = letter;
        controller = ctrl;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        controller.StartSelecting(this);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        controller.HoverSelecting(this);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        controller.FinishSelecting();
    }
}