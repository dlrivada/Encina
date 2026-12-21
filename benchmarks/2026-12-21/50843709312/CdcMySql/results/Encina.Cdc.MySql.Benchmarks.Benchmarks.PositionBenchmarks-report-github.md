```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.82 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |   4.537 ns |  0.2281 ns | 0.0125 ns |  0.66 |    0.01 |      - |         - |        0.00 |
| CreateGtidPosition   |   6.859 ns |  2.6572 ns | 0.1456 ns |  1.00 |    0.00 | 0.0005 |      40 B |        1.00 |
| FromBytes            | 569.820 ns | 75.8571 ns | 4.1580 ns | 83.10 |    1.60 | 0.0076 |     688 B |       17.20 |
| ToBytes              | 656.690 ns | 12.6561 ns | 0.6937 ns | 95.77 |    1.74 | 0.0057 |     504 B |       12.60 |
