```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.04 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean         | Error       | StdDev    | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-------------:|------------:|----------:|-------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |     5.718 ns |   0.9723 ns | 0.0533 ns |   0.75 |    0.01 |      - |         - |        0.00 |
| CreateGtidPosition   |     7.659 ns |   0.8093 ns | 0.0444 ns |   1.00 |    0.00 | 0.0024 |      40 B |        1.00 |
| FromBytes            |   789.616 ns | 173.6523 ns | 9.5185 ns | 103.10 |    1.19 | 0.0410 |     688 B |       17.20 |
| ToBytes              | 1,114.724 ns |  43.8509 ns | 2.4036 ns | 145.54 |    0.78 | 0.0286 |     504 B |       12.60 |
