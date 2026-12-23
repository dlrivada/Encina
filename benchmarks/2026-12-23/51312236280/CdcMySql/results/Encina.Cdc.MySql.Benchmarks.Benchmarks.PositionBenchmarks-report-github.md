```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.98 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean         | Error       | StdDev    | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-------------:|------------:|----------:|-------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |     5.692 ns |   0.5106 ns | 0.0280 ns |   0.74 |    0.00 |      - |         - |        0.00 |
| CreateGtidPosition   |     7.688 ns |   0.1315 ns | 0.0072 ns |   1.00 |    0.00 | 0.0024 |      40 B |        1.00 |
| FromBytes            |   779.606 ns | 136.4443 ns | 7.4790 ns | 101.40 |    0.85 | 0.0410 |     688 B |       17.20 |
| ToBytes              | 1,097.615 ns |  76.1806 ns | 4.1757 ns | 142.77 |    0.48 | 0.0286 |     504 B |       12.60 |
