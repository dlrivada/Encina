```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.64GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.69 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean         | Error       | StdDev    | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-------------:|------------:|----------:|-------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |     5.690 ns |   0.8250 ns | 0.0452 ns |   0.70 |    0.01 |      - |         - |        0.00 |
| CreateGtidPosition   |     8.163 ns |   3.0559 ns | 0.1675 ns |   1.00 |    0.00 | 0.0024 |      40 B |        1.00 |
| FromBytes            |   808.983 ns | 127.2277 ns | 6.9738 ns |  99.13 |    1.90 | 0.0410 |     688 B |       17.20 |
| ToBytes              | 1,088.554 ns |  18.4795 ns | 1.0129 ns | 133.38 |    2.35 | 0.0286 |     504 B |       12.60 |
