```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.43GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.2 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |   4.544 ns |  0.2467 ns | 0.0135 ns |  0.54 |    0.01 |      - |         - |        0.00 |
| CreateGtidPosition   |   8.440 ns |  2.3334 ns | 0.1279 ns |  1.00 |    0.00 | 0.0005 |      40 B |        1.00 |
| FromBytes            | 583.401 ns | 10.8338 ns | 0.5938 ns | 69.13 |    0.91 | 0.0076 |     688 B |       17.20 |
| ToBytes              | 674.143 ns | 40.7114 ns | 2.2315 ns | 79.89 |    1.08 | 0.0057 |     504 B |       12.60 |
