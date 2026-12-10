```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.63GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.46 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean         | Error      | StdDev    | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-------------:|-----------:|----------:|-------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |     5.787 ns |  3.5836 ns | 0.1964 ns |   0.74 |    0.02 |      - |         - |        0.00 |
| CreateGtidPosition   |     7.832 ns |  0.7280 ns | 0.0399 ns |   1.00 |    0.00 | 0.0024 |      40 B |        1.00 |
| FromBytes            |   793.558 ns | 96.3801 ns | 5.2829 ns | 101.32 |    0.73 | 0.0410 |     688 B |       17.20 |
| ToBytes              | 1,062.062 ns | 89.5830 ns | 4.9103 ns | 135.60 |    0.81 | 0.0286 |     504 B |       12.60 |
