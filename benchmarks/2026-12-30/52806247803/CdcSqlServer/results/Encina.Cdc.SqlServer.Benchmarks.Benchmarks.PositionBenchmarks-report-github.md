```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.01GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.63 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| ComparePositions | 3.037 ns | 0.0087 ns | 0.0005 ns |  0.42 |      - |         - |        0.00 |
| CreatePosition   | 7.225 ns | 1.1316 ns | 0.0620 ns |  1.00 | 0.0003 |      24 B |        1.00 |
| FromBytes        | 7.638 ns | 0.6302 ns | 0.0345 ns |  1.06 | 0.0003 |      24 B |        1.00 |
| ToBytes          | 7.271 ns | 0.8499 ns | 0.0466 ns |  1.01 | 0.0004 |      32 B |        1.33 |
