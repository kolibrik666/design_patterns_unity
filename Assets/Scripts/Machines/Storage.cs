using System.Collections.Generic;
using Flyweight;
using UnityEngine;

namespace Machines
{
    public class Storage : Machine
    {
        public override void OnPlaced() 
        {
            base.OnPlaced();
            Debug.Log("Storage placed and ready to receive products.");
        }

        public override void OnRemoved() 
        {
            base.OnRemoved();
        }
        
        /// <summary>
        /// Override to receive products from conveyors and add them to inventory
        /// </summary>
        public override void ReceiveItem(ProductFlyweight productFlyweight) 
        {
            if (productFlyweight == null) 
            {
                Debug.LogWarning("[Storage] Received null product flyweight.");
                return;
            }
            
            var productData = productFlyweight.ProductData;
            
            // Return visual flyweight to pool (storage doesn't need visual representation)
            FlyweightFactory.ReturnToPool(productFlyweight);
            
            if (productData == null) 
            {
                Debug.LogWarning("[Storage] Product flyweight has null ProductData.");
                return;
            }
            
            // Add product to global inventory
            if (InventoryManager.Instance != null) 
            {
                InventoryManager.Instance.AddProduct(productData, 1);
                Debug.Log($"[Storage] Added {productData.ProductName} to inventory.");
            } 
            else 
            {
                Debug.LogError("[Storage] InventoryManager instance not found!");
            }
        }
        
        public override bool CanReceiveItem(ProductData productData) 
        {
            return productData != null && InventoryManager.Instance != null;
        }
    }
}
