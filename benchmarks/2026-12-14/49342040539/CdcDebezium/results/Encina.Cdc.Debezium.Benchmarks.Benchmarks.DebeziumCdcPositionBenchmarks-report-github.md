```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.31GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.43 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method         | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------- |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreatePosition |  4.881 ns |  4.178 ns | 0.2290 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes      | 28.589 ns | 14.810 ns | 0.8118 ns |  5.87 |    0.27 | 0.0181 |     304 B |       12.67 |
| ToBytes        | 22.341 ns | 20.526 ns | 1.1251 ns |  4.58 |    0.27 | 0.0091 |     152 B |        6.33 |
