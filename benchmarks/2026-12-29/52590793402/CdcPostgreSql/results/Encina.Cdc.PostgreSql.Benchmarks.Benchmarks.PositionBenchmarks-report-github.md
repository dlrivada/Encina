```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 0.80GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.69 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| ComparePositions | 2.788 ns | 0.4317 ns | 0.0237 ns |  0.34 |      - |         - |        0.00 |
| CreatePosition   | 8.086 ns | 0.9255 ns | 0.0507 ns |  1.00 | 0.0010 |      24 B |        1.00 |
| FromBytes        | 8.248 ns | 0.5458 ns | 0.0299 ns |  1.02 | 0.0010 |      24 B |        1.00 |
| ToBytes          | 9.873 ns | 1.4994 ns | 0.0822 ns |  1.22 | 0.0013 |      32 B |        1.33 |
