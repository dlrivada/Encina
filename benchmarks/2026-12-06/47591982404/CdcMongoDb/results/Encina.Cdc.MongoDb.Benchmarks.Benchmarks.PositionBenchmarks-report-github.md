```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.82 GB Available
.NET SDK 11.0.100
  [Host]    : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method           | Mean       | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 101.467 ns | 0.4265 ns | 0.6252 ns | 17.68 |    0.27 | 0.0057 |      96 B |        4.00 |
| CreatePosition   |   5.742 ns | 0.0592 ns | 0.0850 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 443.642 ns | 3.2085 ns | 4.7030 ns | 77.28 |    1.36 | 0.0610 |    1024 B |       42.67 |
| ToBytes          | 394.311 ns | 2.6463 ns | 3.7953 ns | 68.69 |    1.17 | 0.0601 |    1008 B |       42.00 |
