```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.96 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean       | Error       | StdDev    | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-----------:|------------:|----------:|-------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |   4.145 ns |   0.4022 ns | 0.0220 ns |   0.54 |    0.00 |      - |         - |        0.00 |
| CreateGtidPosition   |   7.697 ns |   0.4103 ns | 0.0225 ns |   1.00 |    0.00 | 0.0024 |      40 B |        1.00 |
| FromBytes            | 573.625 ns |  77.3353 ns | 4.2390 ns |  74.53 |    0.51 | 0.0410 |     688 B |       17.20 |
| ToBytes              | 790.331 ns | 107.7459 ns | 5.9059 ns | 102.68 |    0.71 | 0.0296 |     504 B |       12.60 |
