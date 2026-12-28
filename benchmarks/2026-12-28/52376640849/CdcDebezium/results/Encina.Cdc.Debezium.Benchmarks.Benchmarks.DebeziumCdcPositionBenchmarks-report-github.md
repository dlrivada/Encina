```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.45 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method         | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------- |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreatePosition |  6.662 ns | 0.5695 ns | 0.0312 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes      | 38.451 ns | 7.7342 ns | 0.4239 ns |  5.77 |    0.06 | 0.0181 |     304 B |       12.67 |
| ToBytes        | 31.008 ns | 3.5813 ns | 0.1963 ns |  4.65 |    0.03 | 0.0091 |     152 B |        6.33 |
