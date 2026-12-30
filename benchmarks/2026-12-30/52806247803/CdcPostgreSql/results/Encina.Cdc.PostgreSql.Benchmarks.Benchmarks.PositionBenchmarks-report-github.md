```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.68 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.502 ns | 0.1789 ns | 0.0098 ns |  0.48 |    0.01 |      - |         - |        0.00 |
| CreatePosition   | 5.244 ns | 2.3306 ns | 0.1277 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 6.508 ns | 0.5721 ns | 0.0314 ns |  1.24 |    0.03 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 7.021 ns | 0.4607 ns | 0.0253 ns |  1.34 |    0.03 | 0.0019 |      32 B |        1.33 |
