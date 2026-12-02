```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.8 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| ComparePositions | 3.179 ns | 0.0824 ns | 0.0045 ns |  0.40 |      - |         - |        0.00 |
| CreatePosition   | 7.984 ns | 0.7331 ns | 0.0402 ns |  1.00 | 0.0003 |      24 B |        1.00 |
| FromBytes        | 9.451 ns | 2.2019 ns | 0.1207 ns |  1.18 | 0.0003 |      24 B |        1.00 |
| ToBytes          | 9.710 ns | 1.0583 ns | 0.0580 ns |  1.22 | 0.0004 |      32 B |        1.33 |
