```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.13 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method           | Mean         | Error      | StdDev     | Median       | Gen0   | Allocated |
|----------------- |-------------:|-----------:|-----------:|-------------:|-------:|----------:|
| ComparePositions |     4.830 ns |  0.0107 ns |  0.0154 ns |     4.826 ns |      - |         - |
| FromBytes        | 2,114.819 ns | 15.2194 ns | 21.8273 ns | 2,117.398 ns | 0.0076 |     744 B |
| ToBytes          |   784.891 ns | 11.5656 ns | 16.2133 ns |   774.704 ns | 0.0029 |     264 B |
