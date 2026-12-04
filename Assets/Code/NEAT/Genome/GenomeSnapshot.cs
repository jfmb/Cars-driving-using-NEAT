using System;
using System.Collections.Generic;

namespace NeatCore.Genetics
{
    [Serializable]
    public sealed class GenomeSnapshot
    {
        public int id;
        public int generation;
        public double fitness;
        public double adjustedFitness;
        public int speciesId;
        public NodeGeneSnapshot[] nodeGenes;
        public ConnectionGeneSnapshot[] connectionGenes;

        public static GenomeSnapshot FromGenome(Genome genome)
        {
            if (genome == null)
            {
                throw new ArgumentNullException(nameof(genome));
            }

            var snapshot = new GenomeSnapshot
            {
                id = genome.Id,
                generation = genome.Generation,
                fitness = genome.Fitness,
                adjustedFitness = genome.AdjustedFitness,
                speciesId = genome.SpeciesId,
                nodeGenes = new NodeGeneSnapshot[genome.NodeGenes.Count],
                connectionGenes = new ConnectionGeneSnapshot[genome.ConnectionGenes.Count]
            };

            for (var i = 0; i < genome.NodeGenes.Count; i++)
            {
                var nodeGene = genome.NodeGenes[i];
                snapshot.nodeGenes[i] = new NodeGeneSnapshot { id = nodeGene.Id, type = nodeGene.Type };
            }

            for (var i = 0; i < genome.ConnectionGenes.Count; i++)
            {
                var connectionGene = genome.ConnectionGenes[i];
                snapshot.connectionGenes[i] = new ConnectionGeneSnapshot
                {
                    innovation = connectionGene.Innovation,
                    inNodeId = connectionGene.InNodeId,
                    outNodeId = connectionGene.OutNodeId,
                    weight = connectionGene.Weight,
                    enabled = connectionGene.Enabled
                };
            }

            return snapshot;
        }

        public Genome ToGenome()
        {
            if (nodeGenes == null || connectionGenes == null)
            {
                throw new InvalidOperationException("Genome snapshot gene arrays must not be null.");
            }

            var genome = new Genome(id)
            {
                Generation = generation,
                Fitness = fitness,
                AdjustedFitness = adjustedFitness,
                SpeciesId = speciesId
            };
            var nodeIds = new HashSet<int>();
            foreach (var nodeGene in nodeGenes)
            {
                if (nodeGene == null || !Enum.IsDefined(typeof(NodeType), nodeGene.type) || !nodeIds.Add(nodeGene.id))
                {
                    throw new InvalidOperationException("Genome snapshot contains an invalid or duplicate node gene.");
                }

                genome.NodeGenes.Add(new NodeGene(nodeGene.id, nodeGene.type));
            }

            var innovations = new HashSet<int>();
            foreach (var connectionGene in connectionGenes)
            {
                if (connectionGene == null || !innovations.Add(connectionGene.innovation) ||
                    !nodeIds.Contains(connectionGene.inNodeId) || !nodeIds.Contains(connectionGene.outNodeId) ||
                    float.IsNaN(connectionGene.weight) || float.IsInfinity(connectionGene.weight))
                {
                    throw new InvalidOperationException(
                        "Genome snapshot contains an invalid connection gene or node reference.");
                }

                genome.ConnectionGenes.Add(new ConnectionGene(
                    connectionGene.innovation,
                    connectionGene.inNodeId,
                    connectionGene.outNodeId,
                    connectionGene.weight,
                    connectionGene.enabled));
            }

            return genome;
        }

        public void ValidateShape(int inputCount, int outputCount)
        {
            if (inputCount <= 0 || outputCount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(inputCount), "Network shape counts must be positive.");
            }

            var genome = ToGenome();
            var actualInputCount = 0;
            var actualOutputCount = 0;
            foreach (var nodeGene in genome.NodeGenes)
            {
                if (nodeGene.Type == NodeType.Input)
                {
                    actualInputCount++;
                }
                else if (nodeGene.Type == NodeType.Output)
                {
                    actualOutputCount++;
                }
            }

            if (actualInputCount != inputCount || actualOutputCount != outputCount)
            {
                throw new InvalidOperationException(
                    $"Genome snapshot has {actualInputCount} inputs and {actualOutputCount} outputs; " +
                    $"expected {inputCount} inputs and {outputCount} outputs.");
            }
        }
    }

    [Serializable]
    public sealed class NodeGeneSnapshot
    {
        public int id;
        public NodeType type;
    }

    [Serializable]
    public sealed class ConnectionGeneSnapshot
    {
        public int innovation;
        public int inNodeId;
        public int outNodeId;
        public float weight;
        public bool enabled;
    }
}
