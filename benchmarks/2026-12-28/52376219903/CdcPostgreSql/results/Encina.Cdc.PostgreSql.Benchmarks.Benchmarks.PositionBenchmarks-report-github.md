```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.72GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.63 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| ComparePositions | 2.889 ns | 0.2394 ns | 0.0131 ns |  0.52 |      - |         - |        0.00 |
| CreatePosition   | 5.585 ns | 0.5444 ns | 0.0298 ns |  1.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 7.240 ns | 1.2823 ns | 0.0703 ns |  1.30 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 7.453 ns | 1.1944 ns | 0.0655 ns |  1.33 | 0.0019 |      32 B |        1.33 |
