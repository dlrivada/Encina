```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.87 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method         | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------- |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreatePosition |  7.692 ns |  3.130 ns | 0.1716 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes      | 50.327 ns | 33.300 ns | 1.8253 ns |  6.55 |    0.24 | 0.0181 |     304 B |       12.67 |
| ToBytes        | 42.172 ns |  9.100 ns | 0.4988 ns |  5.48 |    0.12 | 0.0091 |     152 B |        6.33 |
