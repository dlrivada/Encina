```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.5 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |   4.384 ns |  0.1497 ns | 0.0082 ns |  0.60 |    0.02 |      - |         - |        0.00 |
| CreateGtidPosition   |   7.265 ns |  4.1083 ns | 0.2252 ns |  1.00 |    0.00 | 0.0005 |      40 B |        1.00 |
| FromBytes            | 573.822 ns | 54.7399 ns | 3.0005 ns | 79.03 |    2.18 | 0.0076 |     688 B |       17.20 |
| ToBytes              | 680.483 ns | 73.5319 ns | 4.0305 ns | 93.72 |    2.59 | 0.0057 |     504 B |       12.60 |
