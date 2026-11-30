```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.85 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.494 ns | 0.0211 ns | 0.0012 ns |  0.51 |    0.01 |      - |         - |        0.00 |
| CreatePosition   | 4.889 ns | 2.7443 ns | 0.1504 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 6.686 ns | 0.2216 ns | 0.0121 ns |  1.37 |    0.04 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 5.229 ns | 2.3125 ns | 0.1268 ns |  1.07 |    0.04 | 0.0019 |      32 B |        1.33 |
