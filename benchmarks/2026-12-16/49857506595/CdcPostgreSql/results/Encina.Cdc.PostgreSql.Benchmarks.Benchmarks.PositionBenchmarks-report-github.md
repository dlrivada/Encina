```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.73 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| ComparePositions | 3.119 ns | 0.0361 ns | 0.0020 ns |  0.39 |      - |         - |        0.00 |
| CreatePosition   | 8.009 ns | 1.6900 ns | 0.0926 ns |  1.00 | 0.0003 |      24 B |        1.00 |
| FromBytes        | 8.065 ns | 1.1199 ns | 0.0614 ns |  1.01 | 0.0003 |      24 B |        1.00 |
| ToBytes          | 8.892 ns | 0.3986 ns | 0.0218 ns |  1.11 | 0.0004 |      32 B |        1.33 |
