```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.65 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |   4.558 ns |  0.3789 ns | 0.0208 ns |  0.59 |    0.01 |      - |         - |        0.00 |
| CreateGtidPosition   |   7.692 ns |  2.9225 ns | 0.1602 ns |  1.00 |    0.00 | 0.0005 |      40 B |        1.00 |
| FromBytes            | 581.703 ns | 30.4048 ns | 1.6666 ns | 75.64 |    1.37 | 0.0076 |     688 B |       17.20 |
| ToBytes              | 666.127 ns |  3.6568 ns | 0.2004 ns | 86.62 |    1.56 | 0.0057 |     504 B |       12.60 |
