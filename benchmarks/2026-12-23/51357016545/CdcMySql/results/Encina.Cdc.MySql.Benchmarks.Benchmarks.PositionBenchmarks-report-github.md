```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.96GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.01 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean         | Error       | StdDev    | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-------------:|------------:|----------:|-------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |     5.672 ns |   0.0803 ns | 0.0044 ns |   0.70 |    0.01 |      - |         - |        0.00 |
| CreateGtidPosition   |     8.077 ns |   1.6748 ns | 0.0918 ns |   1.00 |    0.00 | 0.0024 |      40 B |        1.00 |
| FromBytes            |   789.824 ns |  51.8837 ns | 2.8439 ns |  97.79 |    1.01 | 0.0410 |     688 B |       17.20 |
| ToBytes              | 1,121.723 ns | 121.6395 ns | 6.6675 ns | 138.88 |    1.54 | 0.0286 |     504 B |       12.60 |
