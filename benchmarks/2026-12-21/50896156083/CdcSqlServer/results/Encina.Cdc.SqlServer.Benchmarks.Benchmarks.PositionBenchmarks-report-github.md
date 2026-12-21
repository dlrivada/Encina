```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| ComparePositions | 2.864 ns | 0.0901 ns | 0.0049 ns |  0.52 |      - |         - |        0.00 |
| CreatePosition   | 5.535 ns | 0.5922 ns | 0.0325 ns |  1.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 7.077 ns | 0.9065 ns | 0.0497 ns |  1.28 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 6.168 ns | 0.5100 ns | 0.0280 ns |  1.11 | 0.0019 |      32 B |        1.33 |
