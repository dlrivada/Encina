```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.14GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.88 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| ComparePositions | 1.951 ns | 0.0862 ns | 0.0047 ns |  0.49 |      - |         - |        0.00 |
| CreatePosition   | 3.979 ns | 0.6423 ns | 0.0352 ns |  1.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 5.055 ns | 0.8327 ns | 0.0456 ns |  1.27 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 5.001 ns | 0.6460 ns | 0.0354 ns |  1.26 | 0.0019 |      32 B |        1.33 |
