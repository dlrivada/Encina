```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.61GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.82 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean         | Error       | StdDev     | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-------------:|------------:|-----------:|-------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |     5.370 ns |   0.1060 ns |  0.0058 ns |   0.69 |    0.03 |      - |         - |        0.00 |
| CreateGtidPosition   |     7.840 ns |   7.3843 ns |  0.4048 ns |   1.00 |    0.00 | 0.0024 |      40 B |        1.00 |
| FromBytes            |   748.424 ns | 189.7984 ns | 10.4035 ns |  95.62 |    4.36 | 0.0410 |     688 B |       17.20 |
| ToBytes              | 1,102.170 ns | 112.4161 ns |  6.1619 ns | 140.82 |    6.23 | 0.0286 |     504 B |       12.60 |
