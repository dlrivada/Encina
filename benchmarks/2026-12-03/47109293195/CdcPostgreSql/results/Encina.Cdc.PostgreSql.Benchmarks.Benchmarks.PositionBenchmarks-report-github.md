```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.83 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.496 ns | 0.1374 ns | 0.0075 ns |  0.50 |    0.00 |      - |         - |        0.00 |
| CreatePosition   | 4.959 ns | 0.6163 ns | 0.0338 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 6.209 ns | 2.8193 ns | 0.1545 ns |  1.25 |    0.03 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 6.512 ns | 0.6624 ns | 0.0363 ns |  1.31 |    0.01 | 0.0019 |      32 B |        1.33 |
