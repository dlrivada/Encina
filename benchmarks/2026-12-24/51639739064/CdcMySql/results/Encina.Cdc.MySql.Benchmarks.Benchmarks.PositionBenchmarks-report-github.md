```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.47GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean       | Error       | StdDev    | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-----------:|------------:|----------:|-------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |   3.068 ns |   0.6246 ns | 0.0342 ns |   0.63 |    0.01 |      - |         - |        0.00 |
| CreateGtidPosition   |   4.840 ns |   1.7707 ns | 0.0971 ns |   1.00 |    0.00 | 0.0024 |      40 B |        1.00 |
| FromBytes            | 441.102 ns | 180.9203 ns | 9.9169 ns |  91.17 |    2.39 | 0.0410 |     688 B |       17.20 |
| ToBytes              | 587.170 ns | 120.1678 ns | 6.5868 ns | 121.36 |    2.43 | 0.0296 |     504 B |       12.60 |
