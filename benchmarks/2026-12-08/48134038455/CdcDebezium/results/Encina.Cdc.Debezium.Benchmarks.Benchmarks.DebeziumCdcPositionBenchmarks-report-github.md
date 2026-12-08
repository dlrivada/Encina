```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.23 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method         | Mean      | Error    | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------- |----------:|---------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreatePosition |  7.061 ns | 1.123 ns | 0.0616 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes      | 47.665 ns | 6.403 ns | 0.3510 ns |  6.75 |    0.07 | 0.0181 |     304 B |       12.67 |
| ToBytes        | 40.151 ns | 7.222 ns | 0.3958 ns |  5.69 |    0.06 | 0.0091 |     152 B |        6.33 |
