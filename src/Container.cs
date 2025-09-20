namespace ArchLife
{
    public class Container(string name, string type)
    {
        private readonly List<Container> _dependencies = [];

        public string Name { get; } = name;
        public string Type { get; } = type;

        public void AddDependency(Container dependsOn)
        {
            _dependencies.Add(dependsOn);
        }
        public override string ToString()
        {
            return $"{Name}-{Type}: {String.Join(", ", _dependencies.Select(d => d.Name))}";
        }
    }
}
