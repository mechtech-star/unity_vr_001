using UnityEngine;
using UnityEngine.UIElements;

public class MediaPanelController : MonoBehaviour
{
    public UIDocument uiDocument;

    Image mediaImage;
    VisualElement videoContainer;

    void Awake()
    {
        var root = uiDocument.rootVisualElement;
        mediaImage = root.Q<Image>("mediaImage");
        videoContainer = root.Q<VisualElement>("videoContainer");
    }

    public void ShowImage(Texture2D texture)
    {
        videoContainer.AddToClassList("hidden");
        mediaImage.RemoveFromClassList("hidden");

        mediaImage.image = texture;
    }

    public void Hide()
    {
        mediaImage.AddToClassList("hidden");
        videoContainer.AddToClassList("hidden");
    }
}
