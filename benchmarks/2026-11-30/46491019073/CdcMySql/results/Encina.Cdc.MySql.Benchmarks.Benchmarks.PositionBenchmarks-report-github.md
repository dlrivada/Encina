```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.18GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.83 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean         | Error       | StdDev    | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-------------:|------------:|----------:|-------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |     5.683 ns |   0.3294 ns | 0.0181 ns |   0.70 |    0.01 |      - |         - |        0.00 |
| CreateGtidPosition   |     8.177 ns |   1.1554 ns | 0.0633 ns |   1.00 |    0.00 | 0.0024 |      40 B |        1.00 |
| FromBytes            |   762.977 ns | 103.9508 ns | 5.6979 ns |  93.31 |    0.87 | 0.0410 |     688 B |       17.20 |
| ToBytes              | 1,214.658 ns | 119.2716 ns | 6.5377 ns | 148.55 |    1.21 | 0.0286 |     504 B |       12.60 |
