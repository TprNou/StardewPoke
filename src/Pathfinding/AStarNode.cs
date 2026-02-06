using Microsoft.Xna.Framework;

namespace StardewPoke;

public class AStarNode {
  public Point Position { get; }
  public AStarNode Parent { get; set; }
  public int GCost { get; set; }
  public int HCost { get; set; }
  public int FCost => GCost + HCost;
  public AStarNode(Point position, AStarNode parent = null) {
    Position = position;
    Parent = parent;
    GCost = 0;
    HCost = 0;
  }
  public override bool Equals(object obj) {
    return obj is AStarNode other && Position.Equals(other.Position);
  }
  public override int GetHashCode() {
    return Position.GetHashCode();
  }
}
