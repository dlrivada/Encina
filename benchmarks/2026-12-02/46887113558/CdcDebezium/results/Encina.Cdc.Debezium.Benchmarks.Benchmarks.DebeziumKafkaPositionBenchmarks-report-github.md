```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.87GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.68 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean         | Error        | StdDev     | Gen0   | Allocated |
|----------------- |-------------:|-------------:|-----------:|-------:|----------:|
| ComparePositions |     5.443 ns |     2.979 ns |  0.1633 ns |      - |         - |
| FromBytes        | 1,952.249 ns | 1,055.401 ns | 57.8501 ns | 0.0439 |     744 B |
| ToBytes          |   807.597 ns |    25.535 ns |  1.3997 ns | 0.0153 |     264 B |
