```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.56 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.409 ns | 0.0815 ns | 0.0045 ns |  0.46 |    0.00 |      - |         - |        0.00 |
| CreatePosition   | 5.206 ns | 0.0887 ns | 0.0049 ns |  1.00 |    0.00 | 0.0003 |      24 B |        1.00 |
| FromBytes        | 6.242 ns | 2.3017 ns | 0.1262 ns |  1.20 |    0.02 | 0.0003 |      24 B |        1.00 |
| ToBytes          | 5.126 ns | 0.8986 ns | 0.0493 ns |  0.98 |    0.01 | 0.0004 |      32 B |        1.33 |
