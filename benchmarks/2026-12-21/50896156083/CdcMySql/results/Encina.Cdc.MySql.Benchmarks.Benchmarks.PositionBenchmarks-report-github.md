```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.01 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean         | Error       | StdDev    | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-------------:|------------:|----------:|-------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |     5.691 ns |   0.4399 ns | 0.0241 ns |   0.71 |    0.01 |      - |         - |        0.00 |
| CreateGtidPosition   |     7.975 ns |   3.1531 ns | 0.1728 ns |   1.00 |    0.00 | 0.0024 |      40 B |        1.00 |
| FromBytes            |   796.514 ns |  82.3347 ns | 4.5130 ns |  99.91 |    1.93 | 0.0410 |     688 B |       17.20 |
| ToBytes              | 1,151.193 ns | 121.9878 ns | 6.6866 ns | 144.40 |    2.80 | 0.0286 |     504 B |       12.60 |
