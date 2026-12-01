```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.36GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.87 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 1.890 ns | 0.1359 ns | 0.0074 ns |  0.50 |    0.00 |      - |         - |        0.00 |
| CreatePosition   | 3.791 ns | 0.1339 ns | 0.0073 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 4.900 ns | 2.0239 ns | 0.1109 ns |  1.29 |    0.03 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 3.851 ns | 0.2929 ns | 0.0161 ns |  1.02 |    0.00 | 0.0019 |      32 B |        1.33 |
