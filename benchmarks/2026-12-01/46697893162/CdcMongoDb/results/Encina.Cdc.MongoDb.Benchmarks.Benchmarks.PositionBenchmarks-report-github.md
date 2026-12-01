```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.75 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 105.015 ns | 18.722 ns | 1.0262 ns | 16.39 |    0.19 | 0.0057 |      96 B |        4.00 |
| CreatePosition   |   6.407 ns |  1.043 ns | 0.0572 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 440.804 ns | 27.208 ns | 1.4914 ns | 68.81 |    0.57 | 0.0610 |    1024 B |       42.67 |
| ToBytes          | 397.069 ns | 25.742 ns | 1.4110 ns | 61.98 |    0.52 | 0.0601 |    1008 B |       42.00 |
