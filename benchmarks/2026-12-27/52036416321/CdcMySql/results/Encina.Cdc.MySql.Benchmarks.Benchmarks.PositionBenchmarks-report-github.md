```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.08 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method               | Mean         | Error     | StdDev    | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-------------:|----------:|----------:|-------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |     5.674 ns | 0.0145 ns | 0.0203 ns |   0.73 |    0.01 |      - |         - |        0.00 |
| CreateGtidPosition   |     7.827 ns | 0.0768 ns | 0.1026 ns |   1.00 |    0.00 | 0.0024 |      40 B |        1.00 |
| FromBytes            |   780.059 ns | 3.1102 ns | 4.3600 ns |  99.68 |    1.39 | 0.0410 |     688 B |       17.20 |
| ToBytes              | 1,113.854 ns | 5.4296 ns | 7.6115 ns | 142.33 |    2.06 | 0.0286 |     504 B |       12.60 |
