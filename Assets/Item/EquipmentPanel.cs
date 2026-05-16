using System;
using Unity.VisualScripting;
using UnityEngine;

public class EquipmentPanel : MonoBehaviour
{
    [SerializeField] Transform EquipmentSlotParent;
    [SerializeField] EquipmentSlot[] equipmentSlots;

    public event Action<Item> OnItemRightClickedEvent;

    private void Start()
    {
        for (int i = 0; i < equipmentSlots.Length; i ++)
        {
            equipmentSlots[i].OnRightClickEvent += OnItemRightClickedEvent;
        }
    }
    private void OnValidate()
    {
        equipmentSlots = EquipmentSlotParent.GetComponentsInChildren<EquipmentSlot>();  
    }

    public bool AddItem(EquippableItem item, out EquippableItem previousItem)
    {
        for (int i = 0; i < equipmentSlots.Length; i++)
        {
            if (equipmentSlots[i].EquipmentType == item.EquipmentType)
            {
                previousItem = (EquippableItem)equipmentSlots[i].Item;
                equipmentSlots[i].Item = item;
                return true;
            }
            
        }
        previousItem = null;
        return false;
    }



    public bool RemoveItem(EquippableItem item)
    {
        for (int i= 0; i< equipmentSlots.Length; i++)
        {
            if (equipmentSlots[i].EquipmentType == item.EquipmentType)
            {
                equipmentSlots[i].Item = null;
                return true;
            }
        }
        return false;
        
    }
}
