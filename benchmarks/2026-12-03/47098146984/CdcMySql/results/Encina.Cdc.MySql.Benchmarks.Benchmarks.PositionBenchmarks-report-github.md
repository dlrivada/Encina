```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.9 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean       | Error      | StdDev    | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-----------:|-----------:|----------:|-------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |   3.944 ns |  2.0460 ns | 0.1121 ns |   0.61 |    0.02 |      - |         - |        0.00 |
| CreateGtidPosition   |   6.426 ns |  0.6957 ns | 0.0381 ns |   1.00 |    0.00 | 0.0024 |      40 B |        1.00 |
| FromBytes            | 537.899 ns | 21.0480 ns | 1.1537 ns |  83.71 |    0.46 | 0.0410 |     688 B |       17.20 |
| ToBytes              | 798.931 ns | 94.3830 ns | 5.1734 ns | 124.33 |    0.95 | 0.0296 |     504 B |       12.60 |
