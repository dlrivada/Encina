```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.59GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.86 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.525 ns | 1.0591 ns | 0.0581 ns |  0.53 |    0.02 |      - |         - |        0.00 |
| CreatePosition   | 4.805 ns | 2.4400 ns | 0.1337 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 6.087 ns | 1.4082 ns | 0.0772 ns |  1.27 |    0.03 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 7.310 ns | 0.5825 ns | 0.0319 ns |  1.52 |    0.04 | 0.0019 |      32 B |        1.33 |
