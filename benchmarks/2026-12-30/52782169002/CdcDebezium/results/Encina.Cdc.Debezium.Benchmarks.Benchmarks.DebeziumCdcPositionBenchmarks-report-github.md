```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.67GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.37 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method         | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------- |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreatePosition |  6.635 ns | 0.0797 ns | 0.0044 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes      | 39.338 ns | 2.1136 ns | 0.1159 ns |  5.93 |    0.02 | 0.0181 |     304 B |       12.67 |
| ToBytes        | 30.278 ns | 0.6833 ns | 0.0375 ns |  4.56 |    0.01 | 0.0091 |     152 B |        6.33 |
