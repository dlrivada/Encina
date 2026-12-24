```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.88GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.03 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean         | Error       | StdDev    | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-------------:|------------:|----------:|-------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |     5.687 ns |   0.6831 ns | 0.0374 ns |   0.72 |    0.01 |      - |         - |        0.00 |
| CreateGtidPosition   |     7.916 ns |   2.7760 ns | 0.1522 ns |   1.00 |    0.00 | 0.0024 |      40 B |        1.00 |
| FromBytes            |   818.568 ns | 168.4357 ns | 9.2325 ns | 103.43 |    1.99 | 0.0410 |     688 B |       17.20 |
| ToBytes              | 1,088.681 ns |  42.8039 ns | 2.3462 ns | 137.55 |    2.30 | 0.0286 |     504 B |       12.60 |
