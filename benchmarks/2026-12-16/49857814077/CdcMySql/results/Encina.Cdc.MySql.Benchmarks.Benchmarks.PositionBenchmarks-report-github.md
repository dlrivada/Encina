```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.13GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.74 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean         | Error       | StdDev    | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-------------:|------------:|----------:|-------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |     5.664 ns |   0.0457 ns | 0.0025 ns |   0.71 |    0.03 |      - |         - |        0.00 |
| CreateGtidPosition   |     8.002 ns |   6.4110 ns | 0.3514 ns |   1.00 |    0.00 | 0.0024 |      40 B |        1.00 |
| FromBytes            |   800.061 ns |  52.3206 ns | 2.8679 ns | 100.11 |    3.92 | 0.0410 |     688 B |       17.20 |
| ToBytes              | 1,049.699 ns | 128.2672 ns | 7.0308 ns | 131.35 |    5.18 | 0.0286 |     504 B |       12.60 |
