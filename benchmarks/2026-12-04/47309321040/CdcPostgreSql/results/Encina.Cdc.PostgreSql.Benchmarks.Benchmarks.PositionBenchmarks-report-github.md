```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.87 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.501 ns | 0.0841 ns | 0.0046 ns |  0.54 |    0.00 |      - |         - |        0.00 |
| CreatePosition   | 4.664 ns | 0.4932 ns | 0.0270 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 6.071 ns | 1.4572 ns | 0.0799 ns |  1.30 |    0.02 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 6.484 ns | 0.5450 ns | 0.0299 ns |  1.39 |    0.01 | 0.0019 |      32 B |        1.33 |
