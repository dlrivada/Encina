```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.75 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |-----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 102.558 ns |  6.2665 ns | 0.3435 ns | 17.18 |    0.14 | 0.0057 |      96 B |        4.00 |
| CreatePosition   |   5.969 ns |  0.9188 ns | 0.0504 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 466.667 ns | 56.3959 ns | 3.0913 ns | 78.18 |    0.73 | 0.0610 |    1024 B |       42.67 |
| ToBytes          | 428.182 ns | 11.2632 ns | 0.6174 ns | 71.74 |    0.53 | 0.0601 |    1008 B |       42.00 |
