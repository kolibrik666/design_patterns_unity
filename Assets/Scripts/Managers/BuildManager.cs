using System;
using System.Collections.Generic;
using System.Linq;

using Persistence;
using UnityEngine;

using Random = UnityEngine.Random;

public class BuildManager : PersistentSingleton<BuildManager>, IPreSave, IBind<BuildablesStateData>
{
    [field: SerializeField] public SerializableGuid Id { get; set; }
    [SerializeField] private GameData _gameData;

    private BuildablesStateData _buildablesStateData = new();

    private readonly List<BuildableObject> _buildableObjects = new();
    private readonly List<ProductData> _avainableProducts = new();

    public BuildablesStateData BuildablesStateData => _buildablesStateData;

    public List<ProductData> AvainableProducts => _avainableProducts;

    //TODO BuildManager nema mat produkty, tie ma mat Inventory System, BuildManager ma mat iba buildable objekty, ktore maju produkty (Shelf)

    public Transform CanGetProduct(ProductData productData)
    {
        if (productData == null)
        {
            return null;
        }

        CleanupDestroyedBuildables();

        for (int i = 0; i < _buildableObjects.Count; i++)
        {
            if (_buildableObjects[i] is not Shelf shelf || shelf == null)
            {
                continue;
            }

            try
            {
                if (!shelf.CanGetProduct(productData))
                {
                    continue;
                }

                Transform shelfTransform = shelf.transform;
                if (shelfTransform != null)
                {
                    return shelfTransform;
                }
            }
            catch (MissingReferenceException)
            {
                continue;
            }
        }

        return null;
    }

    public bool TryGetProduct(ProductData productData)
    {
        if (productData == null)
        {
            return false;
        }

        CleanupDestroyedBuildables();
        CleanupNullProducts();

        if (!_avainableProducts.Contains(productData))
        {
            return false;
        }

        for (int i = 0; i < _buildableObjects.Count; i++)
        {
            if (_buildableObjects[i] is not Shelf shelf || shelf == null)
            {
                continue;
            }

            try
            {
                if (shelf.TryRemoveProduct(productData))
                {
                    return true;
                }
            }
            catch (MissingReferenceException)
            {
                continue;
            }
        }

        Debug.LogError($"Product {productData.name} not found in available products or shelves.");
        return false;
    }

    public void Bind(BuildablesStateData data)
    {
        var existingBuildables = FindObjectsByType<BuildableObject>(FindObjectsSortMode.None);
        foreach (BuildableObject buildableObject in existingBuildables)
        {
            if (buildableObject != null)
            {
                buildableObject.gameObject.SetActive(false);
                Destroy(buildableObject.gameObject);
            }
        }

        _buildableObjects.Clear();
        _avainableProducts.Clear();
        _buildablesStateData = data ?? CreateEmptyStateData();
        _buildablesStateData.Shelfs ??= new List<ShelfStateData>();
        _buildablesStateData.Buildables ??= new List<BuildableStateData>();

        foreach (BuildableStateData buildableStateData in _buildablesStateData.Buildables)
        {
            if (buildableStateData is ShelfStateData)
            {
                continue;
            }

            TryRestoreBuildable(buildableStateData, out _);
        }

        foreach (ShelfStateData shelf in _buildablesStateData.Shelfs)
        {
            if (!TryRestoreBuildable(shelf, out BuildableObject restoredBuildable))
            {
                continue;
            }

            if (restoredBuildable is not Shelf shelfObject)
            {
                Debug.LogWarning($"Restored buildable is not Shelf for id: {shelf.Id}.");
                GridManager.Instance.RemoveObject(restoredBuildable);
                continue;
            }

            shelf.Sections ??= new List<ShelfSectionStateData>();

            foreach (ShelfSectionStateData sectionData in shelf.Sections)
            {
                ShelfSection section = shelfObject.GetSection(sectionData.Index);
                if (section == null)
                {
                    continue;
                }

                section.Id = sectionData.Id;
                foreach (ProductData product in GetProductsToRestore(sectionData))
                {
                    section.AddProducts(product);
                }
            }
        }

        GridManager.Instance.RebuildNavMesh();
    }

    public void PreSaveData()
    {
        CleanupDestroyedBuildables();

        _buildablesStateData ??= CreateEmptyStateData();
        _buildablesStateData.Shelfs ??= new List<ShelfStateData>();
        _buildablesStateData.Buildables ??= new List<BuildableStateData>();
        _buildablesStateData.Shelfs.Clear();
        _buildablesStateData.Buildables.Clear();

        var uniqueBuildables = _buildableObjects
            .Where(buildable => buildable != null)
            .Distinct();

        foreach (BuildableObject buildableObject in uniqueBuildables)
        {
            if (buildableObject.BuildableData == null)
            {
                Debug.LogWarning($"Skipping save for buildable '{buildableObject.name}' because BuildableData is null.");
                continue;
            }

            if (buildableObject is not Shelf shelf)
            {
                var buildableStateData = new BuildableStateData
                {
                    Id = buildableObject.Id,
                    BuildableData = buildableObject.BuildableData,
                    BuildableDataId = buildableObject.BuildableData.Id,
                    GridPosition = buildableObject.GridPosition,
                    Rotation = buildableObject.Rotation,
                };

                _buildablesStateData.Buildables.Add(buildableStateData);
                continue;
            }

            var shelfData = new ShelfStateData
            {
                Id = shelf.Id,
                BuildableData = shelf.BuildableData,
                BuildableDataId = shelf.BuildableData.Id,
                GridPosition = shelf.GridPosition,
                Rotation = shelf.Rotation,
            };

            foreach (ShelfSection section in shelf.Sections)
            {
                var sectionData = new ShelfSectionStateData
                {
                    Id = section.Id,
                    Index = section.SectionIndex,
                    Products = new List<ProductData>(section.Products.Select(p => p.Item2)),
                    ProductIds = new List<SerializableGuid>(section.Products.Select(p => p.Item2?.FlyweightID ?? SerializableGuid.Empty)),
                };
                shelfData.Sections.Add(sectionData);
            }

            _buildablesStateData.Shelfs.Add(shelfData);
        }
    }

    public bool IsBuildableRegistered(BuildableObject obj)
    {
        CleanupDestroyedBuildables();
        return _buildableObjects.Contains(obj);
    }

    public void RegisterProduct(ProductData productData)
    {
        if (productData == null)
        {
            return;
        }

        if (!_avainableProducts.Contains(productData))
        {
            _avainableProducts.Add(productData);
        }
    }

    public void UnregisterProduct(ProductData productData)
    {
        if (productData == null)
        {
            return;
        }

        _avainableProducts.Remove(productData);
    }

    public void RegisterBuildableObject(BuildableObject obj)
    {
        CleanupDestroyedBuildables();

        if (obj == null || _buildableObjects.Contains(obj))
        {
            return;
        }

        _buildableObjects.Add(obj);
    }

    public void UnregisterBuildableObject(BuildableObject obj)
    {
        if (obj == null)
        {
            return;
        }

        _buildableObjects.Remove(obj);
    }

    public BuildableObject TryGetBuildableById(SerializableGuid id)
    {
        CleanupDestroyedBuildables();

        if (_buildableObjects.Count == 0)
        {
            return null;
        }

        return _buildableObjects.FirstOrDefault(buildable => buildable.Id == id);
    }

    public ProductData TryGetRandomProduct()
    {
        CleanupNullProducts();

        if (_avainableProducts.Count == 0)
        {
            return null;
        }

        int randomIndex = Random.Range(0, _avainableProducts.Count);
        return _avainableProducts[randomIndex];
    }

    private void CleanupDestroyedBuildables()
    {
        for (int i = _buildableObjects.Count - 1; i >= 0; i--)
        {
            if (_buildableObjects[i] != null)
            {
                continue;
            }

            _buildableObjects.RemoveAt(i);
        }
    }

    private BuildablesStateData CreateEmptyStateData()
    {
        return new BuildablesStateData
        {
            Id = Id,
            Shelfs = new List<ShelfStateData>(),
            Buildables = new List<BuildableStateData>(),
        };
    }

    private bool TryRestoreBuildable(BuildableStateData buildableStateData, out BuildableObject restoredBuildable)
    {
        restoredBuildable = null;

        if (buildableStateData == null)
        {
            return false;
        }

        if (buildableStateData.BuildableData == null)
        {
            buildableStateData.BuildableData = ResolveBuildableData(buildableStateData.BuildableDataId);
        }

        if (buildableStateData.BuildableData == null)
        {
            Debug.LogWarning($"Skipping buildable restore for id '{buildableStateData.Id}' because BuildableData is null.");
            return false;
        }

        GameObject buildableGameObject = _gameData.BuildingsFactory.CreateBuilding(
            buildableStateData.BuildableData,
            buildableStateData.GridPosition,
            buildableStateData.Rotation
        );

        if (buildableGameObject == null)
        {
            Debug.LogWarning($"Failed to instantiate buildable for id '{buildableStateData.Id}'.");
            return false;
        }

        restoredBuildable = buildableGameObject.GetComponent<BuildableObject>();
        if (restoredBuildable == null)
        {
            Debug.LogError($"Created object '{buildableGameObject.name}' has no BuildableObject component.");
            Destroy(buildableGameObject);
            return false;
        }

        bool wasPlaced = GridManager.Instance.PlaceObject(
            restoredBuildable,
            buildableStateData.GridPosition,
            buildableStateData.Rotation
        );
        if (!wasPlaced)
        {
            Debug.LogWarning($"Failed to place buildable '{restoredBuildable.name}' at '{buildableStateData.GridPosition}'.");
            Destroy(buildableGameObject);
            restoredBuildable = null;
            return false;
        }

        // OnPlaced creates a new guid, restore persisted id afterwards.
        restoredBuildable.Id = buildableStateData.Id;
        return true;
    }

    private IEnumerable<ProductData> GetProductsToRestore(ShelfSectionStateData sectionData)
    {
        if (sectionData == null)
        {
            yield break;
        }

        if (sectionData.ProductIds != null && sectionData.ProductIds.Count > 0)
        {
            foreach (SerializableGuid productId in sectionData.ProductIds)
            {
                ProductData product = ResolveProductData(productId);
                if (product == null)
                {
                    continue;
                }

                yield return product;
            }

            yield break;
        }

        sectionData.Products ??= new List<ProductData>();
        for (int i = 0; i < sectionData.Products.Count; i++)
        {
            ProductData product = sectionData.Products[i];
            if (product == null)
            {
                continue;
            }

            yield return product;
        }
    }

    private BuildableData ResolveBuildableData(SerializableGuid buildableDataId)
    {
        if (buildableDataId == SerializableGuid.Empty)
        {
            return null;
        }

        if (_gameData == null || _gameData.BuildablesData == null)
        {
            return null;
        }

        return _gameData.BuildablesData.FirstOrDefault(
            buildableData => buildableData != null && buildableData.Id == buildableDataId
        );
    }

    private ProductData ResolveProductData(SerializableGuid productDataId)
    {
        if (productDataId == SerializableGuid.Empty)
        {
            return null;
        }

        if (_gameData == null || _gameData.ProductsData == null)
        {
            return null;
        }

        return _gameData.ProductsData.FirstOrDefault(
            productData => productData != null && productData.FlyweightID == productDataId
        );
    }

    private void CleanupNullProducts()
    {
        for (int i = _avainableProducts.Count - 1; i >= 0; i--)
        {
            if (_avainableProducts[i] != null)
            {
                continue;
            }

            _avainableProducts.RemoveAt(i);
        }
    }
}



