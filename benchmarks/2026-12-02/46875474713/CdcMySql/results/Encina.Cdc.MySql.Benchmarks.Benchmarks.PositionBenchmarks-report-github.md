```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.20GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.78 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean         | Error       | StdDev     | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-------------:|------------:|-----------:|-------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |     5.412 ns |   0.2995 ns |  0.0164 ns |   0.71 |    0.00 |      - |         - |        0.00 |
| CreateGtidPosition   |     7.588 ns |   0.8304 ns |  0.0455 ns |   1.00 |    0.00 | 0.0024 |      40 B |        1.00 |
| FromBytes            |   761.298 ns | 191.5817 ns | 10.5012 ns | 100.33 |    1.31 | 0.0410 |     688 B |       17.20 |
| ToBytes              | 1,097.516 ns |  31.5106 ns |  1.7272 ns | 144.65 |    0.78 | 0.0286 |     504 B |       12.60 |
