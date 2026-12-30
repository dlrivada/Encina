```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.62 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.504 ns | 0.4318 ns | 0.0237 ns |  0.50 |    0.00 |      - |         - |        0.00 |
| CreatePosition   | 5.015 ns | 0.3236 ns | 0.0177 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 6.438 ns | 2.2049 ns | 0.1209 ns |  1.28 |    0.02 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 5.305 ns | 2.7561 ns | 0.1511 ns |  1.06 |    0.03 | 0.0019 |      32 B |        1.33 |
