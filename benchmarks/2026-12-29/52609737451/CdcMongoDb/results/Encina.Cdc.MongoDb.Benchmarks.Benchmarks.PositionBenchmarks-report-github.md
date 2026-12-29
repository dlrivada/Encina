```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.65GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.58 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 101.209 ns |  10.821 ns | 0.5931 ns | 16.43 |    0.30 | 0.0057 |      96 B |        4.00 |
| CreatePosition   |   6.162 ns |   2.340 ns | 0.1283 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 437.076 ns | 110.616 ns | 6.0632 ns | 70.95 |    1.53 | 0.0610 |    1024 B |       42.67 |
| ToBytes          | 399.067 ns |  36.167 ns | 1.9824 ns | 64.78 |    1.19 | 0.0601 |    1008 B |       42.00 |
