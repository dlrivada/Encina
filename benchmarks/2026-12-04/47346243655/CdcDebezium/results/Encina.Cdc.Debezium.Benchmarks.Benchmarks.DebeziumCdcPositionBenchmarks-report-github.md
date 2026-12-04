```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.64 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method         | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------- |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreatePosition |  7.521 ns |  1.146 ns | 0.0628 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes      | 51.907 ns | 32.030 ns | 1.7557 ns |  6.90 |    0.21 | 0.0181 |     304 B |       12.67 |
| ToBytes        | 41.140 ns |  6.719 ns | 0.3683 ns |  5.47 |    0.06 | 0.0091 |     152 B |        6.33 |
