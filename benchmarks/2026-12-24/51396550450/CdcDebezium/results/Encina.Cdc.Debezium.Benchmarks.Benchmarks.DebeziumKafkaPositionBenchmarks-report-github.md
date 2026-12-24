```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.66GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.8 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean         | Error         | StdDev     | Gen0   | Allocated |
|----------------- |-------------:|--------------:|-----------:|-------:|----------:|
| ComparePositions |     5.021 ns |     0.0520 ns |  0.0029 ns |      - |         - |
| FromBytes        | 2,032.103 ns |    26.0842 ns |  1.4298 ns | 0.0420 |     744 B |
| ToBytes          |   932.899 ns | 1,200.0961 ns | 65.7813 ns | 0.0153 |     264 B |
