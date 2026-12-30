```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.23GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.39 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.395 ns | 0.0329 ns | 0.0018 ns |  0.51 |    0.00 |      - |         - |        0.00 |
| CreatePosition   | 4.729 ns | 0.7019 ns | 0.0385 ns |  1.00 |    0.00 | 0.0003 |      24 B |        1.00 |
| FromBytes        | 6.072 ns | 7.0109 ns | 0.3843 ns |  1.28 |    0.07 | 0.0003 |      24 B |        1.00 |
| ToBytes          | 6.469 ns | 6.6308 ns | 0.3635 ns |  1.37 |    0.07 | 0.0004 |      32 B |        1.33 |
