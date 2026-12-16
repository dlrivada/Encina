```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.79GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.74 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 3.228 ns | 0.2237 ns | 0.0123 ns |  0.52 |    0.01 |      - |         - |        0.00 |
| CreatePosition   | 6.170 ns | 2.7285 ns | 0.1496 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 8.573 ns | 1.5547 ns | 0.0852 ns |  1.39 |    0.03 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 8.410 ns | 0.7369 ns | 0.0404 ns |  1.36 |    0.03 | 0.0019 |      32 B |        1.33 |
