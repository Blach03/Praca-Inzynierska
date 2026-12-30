using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class TechNodeUI : MonoBehaviour
{
    public Image backgroundImage;
    public TextMeshProUGUI titleText;
    public Image iconImage;

    private TechnologyNode currentNode;

    public void Setup(TechnologyNode node)
    {
        currentNode = node;

        titleText.text = node.name;

        if (iconImage != null)
        {
            iconImage.enabled = true;
            iconImage.sprite = null;
        }

        if (string.IsNullOrWhiteSpace(node.iconName))
        {
            if (iconImage != null)
            {
                iconImage.enabled = false;
            }
            RefreshColor();
            return;
        }

        ResourceData data = Resources.Load<ResourceData>("Items/" + node.iconName);

        if (data != null)
        {
            if (iconImage != null)
            {
                iconImage.sprite = data.icon;
                iconImage.enabled = data.icon != null;
            }
        }
        else
        {
            Sprite techSprite = Resources.Load<Sprite>("Sprites/" + node.iconName);
            if (techSprite != null)
            {
                if (iconImage != null)
                {
                    iconImage.sprite = techSprite;
                    iconImage.enabled = true;
                }
            }
            else
            {
                if (iconImage != null)
                {
                    iconImage.enabled = false;
                }
            }
        }
        RefreshColor();
    }

    public void RefreshColor()
    {
        if (TechTreeManager.Instance == null) return;

        if (TechTreeManager.Instance.IsResearched(currentNode.id))
        {
            backgroundImage.color = Color.green;
        }
        else if (TechTreeManager.Instance.CanResearch(currentNode))
        {
            backgroundImage.color = new Color(1f, 0.6f, 0f);
        }
        else
        {
            backgroundImage.color = new Color(0.35f, 0.35f, 0.35f, 1f);
        }
    }

    public void OnNodeClicked()
    {
        if (currentNode != null)
        {
            TechDetailsUI.Instance.Open(currentNode);
        }
    }
}
