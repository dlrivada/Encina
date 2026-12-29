```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.03GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.66 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean       | Error      | StdDev    | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-----------:|-----------:|----------:|-------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |   3.229 ns |  0.2723 ns | 0.0149 ns |   0.62 |    0.00 |      - |         - |        0.00 |
| CreateGtidPosition   |   5.177 ns |  0.1770 ns | 0.0097 ns |   1.00 |    0.00 | 0.0024 |      40 B |        1.00 |
| FromBytes            | 457.110 ns | 99.4709 ns | 5.4523 ns |  88.29 |    0.92 | 0.0410 |     688 B |       17.20 |
| ToBytes              | 630.900 ns | 94.3316 ns | 5.1706 ns | 121.86 |    0.89 | 0.0296 |     504 B |       12.60 |
