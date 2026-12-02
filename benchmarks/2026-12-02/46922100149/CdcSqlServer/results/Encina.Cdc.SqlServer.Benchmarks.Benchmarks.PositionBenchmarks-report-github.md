```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.78 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.501 ns | 0.1140 ns | 0.0062 ns |  0.54 |    0.00 |      - |         - |        0.00 |
| CreatePosition   | 4.612 ns | 0.0862 ns | 0.0047 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 6.230 ns | 2.9175 ns | 0.1599 ns |  1.35 |    0.03 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 5.080 ns | 0.6039 ns | 0.0331 ns |  1.10 |    0.01 | 0.0019 |      32 B |        1.33 |
