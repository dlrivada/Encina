```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.62GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.8 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean         | Error       | StdDev     | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-------------:|------------:|-----------:|-------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |     5.682 ns |   0.4886 ns |  0.0268 ns |   0.66 |    0.02 |      - |         - |        0.00 |
| CreateGtidPosition   |     8.659 ns |   4.4685 ns |  0.2449 ns |   1.00 |    0.00 | 0.0024 |      40 B |        1.00 |
| FromBytes            |   784.749 ns | 114.2524 ns |  6.2626 ns |  90.67 |    2.28 | 0.0410 |     688 B |       17.20 |
| ToBytes              | 1,191.548 ns | 206.7104 ns | 11.3305 ns | 137.68 |    3.52 | 0.0286 |     504 B |       12.60 |
