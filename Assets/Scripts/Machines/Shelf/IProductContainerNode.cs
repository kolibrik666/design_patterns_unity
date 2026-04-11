using System.Collections.Generic;

public interface IProductContainerNode
{
    SerializableGuid Id { get; }
    IReadOnlyList<IProductContainerNode> Children { get; }

    bool CanAddProduct(ProductData productData, int quantity);
    bool TryAddProduct(ProductData productData, int quantity, out SerializableGuid targetLeafId);

    bool CanRemoveProduct(ProductData productData, int quantity);
    bool TryRemoveProduct(ProductData productData, int quantity, SerializableGuid preferredLeafId = default);

    int CountProduct(ProductData productData);

    void AddChild(IProductContainerNode child);
    void RemoveChild(IProductContainerNode child);
}