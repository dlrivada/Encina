```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.10GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.64 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| ComparePositions | 3.036 ns | 0.0688 ns | 0.0038 ns |  0.38 |      - |         - |        0.00 |
| CreatePosition   | 7.955 ns | 0.3479 ns | 0.0191 ns |  1.00 | 0.0003 |      24 B |        1.00 |
| FromBytes        | 8.064 ns | 0.4098 ns | 0.0225 ns |  1.01 | 0.0003 |      24 B |        1.00 |
| ToBytes          | 9.964 ns | 1.3016 ns | 0.0713 ns |  1.25 | 0.0004 |      32 B |        1.33 |
