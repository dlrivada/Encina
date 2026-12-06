```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.66 GB Available
.NET SDK 11.0.100
  [Host]    : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method           | Mean         | Error     | StdDev     | Gen0   | Allocated |
|----------------- |-------------:|----------:|-----------:|-------:|----------:|
| ComparePositions |     5.080 ns | 0.0587 ns |  0.0860 ns |      - |         - |
| FromBytes        | 2,048.779 ns | 7.9664 ns | 11.6771 ns | 0.0076 |     744 B |
| ToBytes          |   742.939 ns | 3.9430 ns |  5.7796 ns | 0.0029 |     264 B |
