```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.86GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.82 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 3.217 ns | 0.1545 ns | 0.0085 ns |  0.54 |    0.00 |      - |         - |        0.00 |
| CreatePosition   | 5.964 ns | 0.0391 ns | 0.0021 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 8.017 ns | 4.2153 ns | 0.2311 ns |  1.34 |    0.03 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 7.389 ns | 2.5889 ns | 0.1419 ns |  1.24 |    0.02 | 0.0019 |      32 B |        1.33 |
