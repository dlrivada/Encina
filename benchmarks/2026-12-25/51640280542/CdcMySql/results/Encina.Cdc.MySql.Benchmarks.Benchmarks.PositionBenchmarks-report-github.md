```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.72 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean       | Error       | StdDev     | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-----------:|------------:|-----------:|-------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |   3.011 ns |   0.4495 ns |  0.0246 ns |   0.59 |    0.01 |      - |         - |        0.00 |
| CreateGtidPosition   |   5.092 ns |   1.9043 ns |  0.1044 ns |   1.00 |    0.00 | 0.0024 |      40 B |        1.00 |
| FromBytes            | 438.697 ns | 312.3693 ns | 17.1220 ns |  86.17 |    3.28 | 0.0410 |     688 B |       17.20 |
| ToBytes              | 616.729 ns | 131.6277 ns |  7.2150 ns | 121.15 |    2.46 | 0.0296 |     504 B |       12.60 |
