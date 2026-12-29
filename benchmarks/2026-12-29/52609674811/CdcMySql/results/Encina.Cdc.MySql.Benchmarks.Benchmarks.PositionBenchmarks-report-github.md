```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.7 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean       | Error       | StdDev    | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-----------:|------------:|----------:|-------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |   4.135 ns |   0.0869 ns | 0.0048 ns |   0.63 |    0.00 |      - |         - |        0.00 |
| CreateGtidPosition   |   6.611 ns |   0.1390 ns | 0.0076 ns |   1.00 |    0.00 | 0.0024 |      40 B |        1.00 |
| FromBytes            | 558.079 ns | 156.5907 ns | 8.5833 ns |  84.42 |    1.13 | 0.0410 |     688 B |       17.20 |
| ToBytes              | 776.695 ns |  23.1191 ns | 1.2672 ns | 117.49 |    0.20 | 0.0296 |     504 B |       12.60 |
