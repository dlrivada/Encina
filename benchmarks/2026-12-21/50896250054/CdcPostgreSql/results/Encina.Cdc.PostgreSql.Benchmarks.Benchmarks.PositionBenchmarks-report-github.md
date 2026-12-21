```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.05 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 3.238 ns | 0.6243 ns | 0.0342 ns |  0.54 |    0.01 |      - |         - |        0.00 |
| CreatePosition   | 6.051 ns | 0.7220 ns | 0.0396 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 8.481 ns | 3.1403 ns | 0.1721 ns |  1.40 |    0.03 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 9.036 ns | 1.2340 ns | 0.0676 ns |  1.49 |    0.01 | 0.0019 |      32 B |        1.33 |
