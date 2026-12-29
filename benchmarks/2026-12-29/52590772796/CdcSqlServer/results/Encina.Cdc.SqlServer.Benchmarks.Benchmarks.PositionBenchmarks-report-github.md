```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.65 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.504 ns | 0.1749 ns | 0.0096 ns |  0.52 |    0.01 |      - |         - |        0.00 |
| CreatePosition   | 4.773 ns | 2.7340 ns | 0.1499 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 6.474 ns | 0.9525 ns | 0.0522 ns |  1.36 |    0.04 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 5.087 ns | 0.6037 ns | 0.0331 ns |  1.07 |    0.03 | 0.0019 |      32 B |        1.33 |
